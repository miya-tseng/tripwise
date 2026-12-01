Feature: Plan a new trip with AI
  As a traveler
  I want to tell the AI where and when I want to go
  So that it creates the trip and its itinerary without filling in forms first

  Background:
    Given I counted the trips

  Scenario: The planner proposes a new trip with activities from one sentence
    When I ask the trip planner "2026-12-10 去京都玩 2 天，幫我排行程"
    Then the response status is 200
    And the planner proposes the trip "Kyoto" to "fake-city-kyoto" from 2026-12-10 to 2026-12-11
    And the planner proposes "Add Fushimi Inari Taisha 2026-12-10 09:00-10:30, Add Kiyomizu-dera 2026-12-10 11:00-12:30"
    And the planner replies "我提議了 2 項變更，確認後按下方按鈕套用。"
    And no trip was created

  Scenario: Creating the proposed trip
    Given I asked the trip planner "2026-12-10 去京都玩 2 天"
    When I create the proposed trip
    Then the response status is 201
    And the created trip "Kyoto" is from 2026-12-10 to 2026-12-11 in "Kyoto"
    And the created trip has the activities "Fushimi Inari Taisha, Kiyomizu-dera"

  Scenario: Follow-up messages edit the proposed trip
    Given I asked the trip planner "2026-12-10 去京都玩 2 天"
    When I ask the trip planner "刪除清水寺"
    Then the response status is 200
    And the planner proposes the trip "Kyoto" to "fake-city-kyoto" from 2026-12-10 to 2026-12-11
    And the planner proposes "Add Fushimi Inari Taisha 2026-12-10 09:00-10:30"

  Scenario: The planner asks where when no destination is given
    When I ask the trip planner "想出去玩"
    Then the response status is 200
    And the planner replies "想去哪裡玩呢？告訴我城市和日期，例如「12 月 10 日去京都玩 4 天」。"
    And the planner proposes no trip

  Scenario: The planner replies in English to English
    When I ask the trip planner "Kyoto for 2 days from 2026-12-10"
    Then the response status is 200
    And the planner proposes the trip "Kyoto" to "fake-city-kyoto" from 2026-12-10 to 2026-12-11
    And the planner replies "I proposed 2 changes. Review them and press Apply."

  Scenario: Asking about my trips on the all trips page
    Given a trip "Lisbon" from 2026-06-01 to 2026-06-03 exists
    When I ask the trip planner "How many trips do I have?" on the "Trips" page
    Then the response status is 200
    And the planner replies "This page lists your trips. Tell me where and when you want to go and I will plan a new trip."
    And the planner was told "- Lisbon, 2026-06-01 to 2026-06-03 (3 days)"

  Scenario: A proposed trip that breaks the rules is not created
    When I create a planned trip "Too long" from 2026-12-01 to 2027-02-01
    Then the response status is 400
    And no trip was created
