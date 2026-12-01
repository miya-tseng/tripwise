Feature: Find the places of activities
  As a traveler
  I want activities written by name to be linked to real places
  So that maps, travel times and nearby ideas work for them

  Background:
    Given a trip "Tokyo" from 2021-05-01 to 2021-05-03 exists

  Scenario: Activities without a place are linked by their name
    Given the trip has a Sightseeing activity "Visit Senso-ji" without a place on 2021-05-01 from 09:00 to 10:00
    And the trip has a Food activity "Lunch: Tokyo Skytree" without a place on 2021-05-01 from 12:00 to 13:00
    When I find the places of the activities
    Then the response status is 200
    And the activities "Lunch: Tokyo Skytree" are linked to "Tokyo Skytree"
    And "Visit Senso-ji" could not be found

  Scenario: Activities that are not places are left alone
    Given the trip has an activity "Free time" on 2021-05-01 from 15:00 to 16:00
    When I find the places of the activities
    Then the response status is 200
    And no activity was linked
