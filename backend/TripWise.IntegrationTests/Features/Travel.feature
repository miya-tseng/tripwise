Feature: Travel between places
  As a traveler
  I want to see how to get between consecutive places with distance and travel time
  So that I know whether my day is realistic

  Background:
    Given a trip "Tokyo" from 2021-05-01 to 2021-05-03 exists

  Scenario: Consecutive places show how long it takes to get there
    Given the trip has the place "fake-senso-ji" on 2021-05-01 from 09:00 to 10:00
    And the trip has the place "fake-tokyo-skytree" on 2021-05-01 from 10:30 to 12:00
    When I get the travel between places
    Then the response status is 200
    And the travel is "Senso-ji → Tokyo Skytree: Transit 12 min, 1783 m, gap 30 min"

  Scenario: A connection that is too tight is flagged
    Given the trip has the place "fake-senso-ji" on 2021-05-01 from 09:00 to 10:00
    And the trip has the place "fake-tokyo-skytree" on 2021-05-01 from 10:05 to 12:00
    When I get the travel between places
    Then the travel is "Senso-ji → Tokyo Skytree: Transit 12 min, 1783 m, gap 5 min, not enough time"

  Scenario: Activities without a place are skipped and days are kept apart
    Given the trip has the place "fake-senso-ji" on 2021-05-01 from 09:00 to 10:00
    And the trip has an activity "Lunch" on 2021-05-01 from 12:00 to 13:00
    And the trip has the place "fake-tokyo-skytree" on 2021-05-01 from 14:00 to 15:00
    And the trip has the place "fake-ueno-park" on 2021-05-02 from 09:00 to 10:00
    When I get the travel between places
    Then the travel is "Senso-ji → Tokyo Skytree: Transit 12 min, 1783 m, gap 240 min"

  Scenario: Choosing how to get to a place
    Given the trip has the place "fake-senso-ji" on 2021-05-01 from 09:00 to 10:00
    And the trip has the place "fake-tokyo-skytree" on 2021-05-01 from 10:30 to 12:00
    When I choose to get to "Tokyo Skytree" by "Walk"
    Then the response status is 204
    And the travel is "Senso-ji → Tokyo Skytree: Walk (chosen) 23 min, 1783 m, gap 30 min"

  Scenario: Going back to the trip's default way to travel
    Given the trip has the place "fake-senso-ji" on 2021-05-01 from 09:00 to 10:00
    And the trip has the place "fake-tokyo-skytree" on 2021-05-01 from 10:30 to 12:00
    And I chose to get to "Tokyo Skytree" by "Drive"
    When I choose to get to "Tokyo Skytree" by default
    Then the travel is "Senso-ji → Tokyo Skytree: Transit 12 min, 1783 m, gap 30 min"

  Scenario: Walking is shown for a short way when there is no public transport
    Given the trip has the place "fake-senso-ji" on 2021-05-01 from 09:00 to 10:00
    And the trip has the place "fake-tokyo-skytree" on 2021-05-01 from 10:30 to 12:00
    And public transport routes are not available
    When I get the travel between places
    Then the travel is "Senso-ji → Tokyo Skytree: Walk 23 min, 1783 m, gap 30 min"

  Scenario: Driving is shown for a long way when there is no public transport
    Given the trip has the place "fake-senso-ji" on 2021-05-01 from 09:00 to 10:00
    And the trip has the place "fake-tokyo-tower" on 2021-05-01 from 11:00 to 12:00
    And public transport routes are not available
    When I get the travel between places
    Then the travel is "Senso-ji → Tokyo Tower: Drive 28 min, 10106 m, gap 60 min"

  Scenario: The day starts and ends at the hotel
    Given the trip has a stay at the place "fake-tokyo-tower" from 2021-05-01 to 2021-05-03
    And the trip has the place "fake-senso-ji" on 2021-05-02 from 09:00 to 10:00
    And the trip has the place "fake-tokyo-skytree" on 2021-05-02 from 10:30 to 12:00
    When I get the travel between places
    Then the travel is "Tokyo Tower → Senso-ji: Transit 40 min, 10106 m, gap 0 min | Senso-ji → Tokyo Skytree: Transit 12 min, 1783 m, gap 30 min | Tokyo Skytree → Tokyo Tower: Transit 42 min, 10682 m, gap 0 min"

  Scenario: Choosing how to get to an unknown activity
    When I choose to get to an unknown activity by "Walk"
    Then the response status is 404

  Scenario: Travel for an unknown trip
    When I get the travel of an unknown trip
    Then the response status is 404
