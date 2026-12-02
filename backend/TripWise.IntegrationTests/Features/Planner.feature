Feature: Plan with AI
  As a traveler
  I want to tell an AI agent what trip I want
  So that it builds the itinerary for me

  Background:
    Given a trip "Tokyo" from 2021-05-01 to 2021-05-03 exists
    And the trip has an activity "Breakfast" on 2021-05-01 from 08:00 to 09:00

  Scenario: The planner proposes real places without changing the trip
    When I ask the planner "Add Senso-ji and Tokyo Skytree on day 1"
    Then the response status is 200
    And the planner replies "I proposed 2 changes. Review them and press Apply."
    And the planner proposes "Add Senso-ji 2021-05-01 09:30-11:00, Add Tokyo Skytree 2021-05-01 11:30-13:00"
    And the proposed "Senso-ji" is the real place "fake-senso-ji"
    And the trip has only the activities "Breakfast"

  Scenario: Applying the proposal adds the activities with their places
    Given I asked the planner "Add Senso-ji on day 2"
    When I apply the proposal
    Then the response status is 204
    And the trip has only the activities "Breakfast, Senso-ji"
    And the activity "Senso-ji" is on 2021-05-02 from 09:00 to 10:30 at the place "fake-senso-ji"

  Scenario: The planner is told when there is not enough time to get to the next place
    Given the trip has the place "fake-tokyo-tower" on 2021-05-01 from 09:30 to 11:00
    When I ask the planner "Add Senso-ji on day 1"
    Then the response status is 200
    And the planner proposes "Add Senso-ji 2021-05-01 11:30-13:00"
    And a planner tool said "Travel from Tokyo Tower: 40 min by transit, but only 30 min between them, not enough time."
    And the planner was told "| Senso-ji* | NOT ENOUGH TIME from Tokyo Tower: 40 min by transit, 30 min gap"

  Scenario: The planner moves an activity
    Given I asked the planner "Move Breakfast to day 2 at 08:30"
    When I apply the proposal
    Then the response status is 204
    And the activity "Breakfast" is on 2021-05-02 from 08:30 to 09:30

  Scenario: The planner removes an activity
    Given I asked the planner "Remove Breakfast"
    When I apply the proposal
    Then the response status is 204
    And the trip has no activities

  Scenario: Follow-up messages build on the earlier proposal
    Given I asked the planner "Add Senso-ji on day 1"
    When I ask the planner "Add Tokyo Skytree on day 1"
    Then the response status is 200
    And the planner proposes "Add Senso-ji 2021-05-01 09:30-11:00, Add Tokyo Skytree 2021-05-01 11:30-13:00"
    And the planner was given the conversation "User: Add Senso-ji on day 1 | Assistant: I proposed 1 change. Review them and press Apply. | User: Add Tokyo Skytree on day 1"

  Scenario: The planner understands Chinese and replies in Chinese
    When I ask the planner "把淺草寺加到第 2 天"
    Then the response status is 200
    And the planner proposes "Add Senso-ji 2021-05-02 09:00-10:30"
    And the planner replies "我提議了 1 項變更，確認後按下方按鈕套用。"

  Scenario: Taking back a proposed activity
    Given I asked the planner "Add Senso-ji on day 1"
    When I ask the planner "Remove Senso-ji"
    Then the response status is 200
    And the planner proposes nothing

  Scenario: The planner explains a change that breaks the rules
    When I ask the planner "Move Breakfast to day 9"
    Then the response status is 200
    And the planner replies "I could not change the plan: Activity date must be within the trip dates."
    And the planner proposes nothing

  Scenario: A proposal that breaks the rules is not applied
    When I apply an activity "Coffee" on 2021-05-01 from 08:30 to 09:30
    Then the response status is 409
    And the trip has only the activities "Breakfast"

  Scenario: An empty message is rejected
    When I ask the planner " "
    Then the response status is 400

  Scenario: The planner is unavailable
    Given the planner is unavailable
    When I ask the planner "Add Senso-ji"
    Then the response status is 502
    And the error code is "plannerUnavailable"

  Scenario: Planning an unknown trip
    When I ask the planner about an unknown trip
    Then the response status is 404

  Scenario: Asking what the overview chart means
    Given the trip has an activity "Lunch" on 2021-05-02 from 12:00 to 13:00 costing 500
    When I ask the planner "What does this chart mean?" on the "Overview" page
    Then the response status is 200
    And the planner replies "This page shows where the money goes. The tiles sum up the trip, the spend by day chart stacks activities (blue) and the stay (orange) for each day, and the other cards break the spend down by category, by currency and by the biggest expenses."
    And the planner proposes nothing
    And the planner was told "Spend by day: a stacked bar chart"
    And the planner was told "Total NT$500"
    And the planner was told "Day 2 (2021-05-02) activities NT$500"

  Scenario: Asking about the checklist in Chinese
    When I ask the planner "這頁是什麼意思？" on the "Checklist" page
    Then the response status is 200
    And the planner replies "這頁是待辦清單：上面是行程裡還要訂的活動和住宿，下面是你自己加的要帶、要做的事，做完就打勾。"
    And the planner was told "The checklist page"

  Scenario: Sending too many messages in a minute is limited
    When I ask the planner "Hi" 11 times
    Then the response status is 429
    And the error detail is "That was too many tries in a short time. Please wait a little and try again."
    And the error code is "tooManyRequests"

  Scenario: The planner stops for the day when the daily limit is reached
    Given the planner can make 0 more model calls today
    When I ask the planner "Add Senso-ji on day 1"
    Then the response status is 429
    And the error detail is "The AI planner has reached today's limit. Please try again tomorrow."
    And the error code is "plannerLimitReached"

  Scenario: The planner returns its draft when the daily limit runs out mid-plan
    Given the planner can make 1 more model calls today
    When I ask the planner "Add Senso-ji on day 1"
    Then the response status is 200
    And the planner proposes "Add Senso-ji 2021-05-01 09:30-11:00"
